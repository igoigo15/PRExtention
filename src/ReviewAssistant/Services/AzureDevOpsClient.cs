using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ReviewAssistant.Models;

namespace ReviewAssistant.Services
{
    public class AzureDevOpsClient
    {
        private HttpClient _http;
        private string _organization;
        private string _project;
        private string _repository;
        private string _pat;

        public AzureDevOpsClient()
        {
            _http = new HttpClient();
        }

        public async Task LoadSettingsAsync(Settings.ExtensionSettings settings)
        {
            _organization = settings.Organization;
            _project = settings.Project;
            _repository = settings.Repository;
            _pat = settings.PAT;
            var auth = Convert.ToBase64String(Encoding.ASCII.GetBytes($":{_pat}"));
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            await Task.CompletedTask;
        }

        public static async Task<Settings.ExtensionSettings> LoadSettingsAsync()
        {
            return await Settings.ExtensionSettings.LoadAsync();
        }

        public async Task<Side> DetectSideForFileAsync(string filePath, int pullRequestId)
        {
            try
            {
                var repoId = await GetRepositoryIdAsync(_repository);
                if (string.IsNullOrEmpty(repoId)) return Side.None;

                // Get iterations
                var itersUrl = $"https://dev.azure.com/{_organization}/{_project}/_apis/git/repositories/{repoId}/pullRequests/{pullRequestId}/iterations?api-version=6.0";
                var itersResp = await _http.GetAsync(itersUrl);
                if (!itersResp.IsSuccessStatusCode) return Side.None;
                var itersText = await itersResp.Content.ReadAsStringAsync();
                var itersDoc = JObject.Parse(itersText);
                int latestId = -1;
                if (itersDoc.TryGetValue("value", out var arr))
                {
                    foreach (var v in arr as JArray)
                    {
                        var idToken = v["id"];
                        if (idToken != null && int.TryParse(idToken.ToString(), out int idVal))
                        {
                            if (idVal > latestId) latestId = idVal;
                        }
                    }
                }
                if (latestId < 0) return Side.None;

                // Get changes for latest iteration
                var changesUrl = $"https://dev.azure.com/{_organization}/{_project}/_apis/git/repositories/{repoId}/pullRequests/{pullRequestId}/iterations/{latestId}/changes?api-version=6.0";
                var changesResp = await _http.GetAsync(changesUrl);
                if (!changesResp.IsSuccessStatusCode) return Side.None;
                var changesText = await changesResp.Content.ReadAsStringAsync();
                var changesDoc = JObject.Parse(changesText);

                if (changesDoc.TryGetValue("changes", out var changesArr))
                {
                    foreach (var ch in changesArr as JArray)
                    {
                        var item = ch["item"];
                        var pathEl = item?["path"];
                        if (pathEl != null)
                        {
                            var path = pathEl.ToString();
                            if (string.Equals(NormalizePath(path), NormalizePath(filePath), StringComparison.OrdinalIgnoreCase))
                            {
                                var changeTypeEl = ch["changeType"];
                                var ct = changeTypeEl?.ToString();
                                if (ct != null && ct.IndexOf("delete", StringComparison.OrdinalIgnoreCase) >= 0)
                                    return Side.Left;
                                else
                                    return Side.Right;
                            }
                        }
                    }
                }

                return Side.None;
            }
            catch
            {
                return Side.None;
            }
        }

        private static string NormalizePath(string p)
        {
            if (string.IsNullOrEmpty(p)) return p;
            return p.Replace("\\", "/");
        }

        private async Task<string> GetRepositoryIdAsync(string repositoryName)
        {
            var url = $"https://dev.azure.com/{_organization}/{_project}/_apis/git/repositories/{Uri.EscapeDataString(repositoryName)}?api-version=6.0";
            var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            var text = await resp.Content.ReadAsStringAsync();
            var doc = JObject.Parse(text);
            var idEl = doc["id"];
            if (idEl != null) return idEl.ToString();
            return null;
        }

        public async Task<bool> PostReviewThreadAsync(string project, string repositoryName, int pullRequestId, ReviewItem item)
        {
            var repoId = await GetRepositoryIdAsync(repositoryName);
            if (string.IsNullOrEmpty(repoId)) throw new InvalidOperationException("Repository not found");

            string bodyText;
            var commentText = string.IsNullOrWhiteSpace(item.MyComment) ? item.CopilotFinding : $"{item.CopilotFinding}\n\n{item.MyComment}";

            if (item.Side == Side.None)
            {
                bodyText = $"(参考) 指摘位置: {item.FilePath} L{item.Line}\n\n{commentText}";
                // file comment (no threadContext)
                var postObj = new
                {
                    comments = new[] { new { parentCommentId = 0, content = bodyText, commentType = 1 } }
                };
                var json = JsonConvert.SerializeObject(postObj);
                var url = $"https://dev.azure.com/{_organization}/{project}/_apis/git/repositories/{repoId}/pullRequests/{pullRequestId}/threads?api-version=6.0";
                var resp = await _http.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));
                return resp.IsSuccessStatusCode;
            }
            else
            {
                // line comment using threadContext
                var threadContext = new Dictionary<string, object>
                {
                    ["filePath"] = item.FilePath
                };
                if (item.Side == Side.Right)
                {
                    threadContext["rightFileStart"] = new { line = item.Line, offset = 1 };
                    threadContext["rightFileEnd"] = new { line = item.Line, offset = 1 };
                }
                else
                {
                    threadContext["leftFileStart"] = new { line = item.Line, offset = 1 };
                    threadContext["leftFileEnd"] = new { line = item.Line, offset = 1 };
                }

                var postObj = new
                {
                    comments = new[] { new { parentCommentId = 0, content = commentText, commentType = 1 } },
                    threadContext
                };
                var json = JsonConvert.SerializeObject(postObj);
                var url = $"https://dev.azure.com/{_organization}/{project}/_apis/git/repositories/{repoId}/pullRequests/{pullRequestId}/threads?api-version=6.0";
                var resp = await _http.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));
                return resp.IsSuccessStatusCode;
            }
        }
    }
}