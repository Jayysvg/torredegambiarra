using System;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

namespace TorreDeGambiarra
{
    internal sealed class RankingApi
    {
        [Serializable]
        private sealed class Config
        {
            public string url;
            public string publishableKey;
        }

        [Serializable]
        internal sealed class Entry
        {
            public string nickname;
            public long score;
            public int height;
            public int pieces;
            public bool legacy;
        }

        [Serializable]
        private sealed class Response
        {
            public Entry[] entries;
        }

        [Serializable]
        private sealed class ApiError
        {
            public string code;
        }

        [Serializable]
        internal sealed class Submission
        {
            public string p_run;
            public string p_name;
            public int p_height;
            public int p_pieces;
        }

        private readonly Config config;

        public RankingApi()
        {
            TextAsset asset = Resources.Load<TextAsset>("Ranking");
            config = asset == null ? null : JsonUtility.FromJson<Config>(asset.text);
        }

        public bool Ready => config != null && !string.IsNullOrWhiteSpace(config.url)
            && Uri.TryCreate(config.url.Trim(), UriKind.Absolute, out Uri endpoint)
            && endpoint.Scheme == Uri.UriSchemeHttps && endpoint.AbsolutePath == "/"
            && endpoint.Query.Length == 0 && endpoint.Fragment.Length == 0
            && !string.IsNullOrWhiteSpace(config.publishableKey)
            && config.publishableKey.Trim().StartsWith("sb_publishable_", StringComparison.Ordinal);

        public static bool ValidNickname(string name)
        {
            return Regex.IsMatch(name, @"\A[A-Za-z0-9][A-Za-z0-9 _-]{1,15}\z");
        }

        public IEnumerator Send(Submission submission, Action<Entry[], string> complete, bool legacy = false)
        {
            if (!Ready)
            {
                complete(null, "Ranking online ainda sem configuração.");
                yield break;
            }

            string method = submission == null ? "gambiarra_top" : "gambiarra_submit";
            if (!legacy)
                method += "_v2";
            string endpoint = config.url.Trim().TrimEnd('/') + "/rest/v1/rpc/" + method;
            string body = submission == null ? "{}" : JsonUtility.ToJson(submission);
            using (var request = new UnityWebRequest(endpoint, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("apikey", config.publishableKey.Trim());
                request.timeout = 10;
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    string code = ErrorCode(request.downloadHandler.text);
                    if (!legacy && submission == null && code == "PGRST202")
                    {
                        yield return Send(null, complete, true);
                        yield break;
                    }

                    string message = code == "PGRST202" ? "O ranking ainda precisa da atualização do banco."
                        : code == "22023" || code == "23514" ? "O banco recusou os dados da partida."
                        : "Ranking indisponível. Tente atualizar.";
                    complete(null, message);
                    yield break;
                }

                Response response = null;
                try
                {
                    response = JsonUtility.FromJson<Response>("{\"entries\":" + request.downloadHandler.text + "}");
                }
                catch (ArgumentException)
                {
                    // An unexpected response is handled as a recoverable ranking failure.
                }
                if (legacy && response?.entries != null)
                {
                    foreach (Entry entry in response.entries)
                    {
                        entry.height = (int)entry.score;
                        entry.legacy = true;
                    }
                }
                complete(response?.entries, response?.entries == null ? "Resposta inválida do ranking." : null);
            }
        }
        private static string ErrorCode(string body)
        {
            if (string.IsNullOrEmpty(body))
                return null;
            try
            {
                return JsonUtility.FromJson<ApiError>(body)?.code;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}

