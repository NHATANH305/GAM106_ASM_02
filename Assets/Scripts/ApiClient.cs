using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Collections.Generic;

// DTO map 1-1 với JSON camelCase của GameBackendAPI.
[Serializable] public class LoginRequest { public string username; public string password; }
[Serializable] public class LoginResponse { public string token; public string username; public string role; }
[Serializable] public class AccountDto { public int id; public string username; public string role; public string accountCode; public double balance; }
[Serializable] public class CharacterClassDto { public int id; public string name; public int baseHp; public int baseAttack; public int baseDefense; public int hpPerLevel; public int attackPerLevel; public int defensePerLevel; }
[Serializable] public class CharacterDto { public int id; public string name; public int classId; public string className; public int level; public int hp; public int attack; public int defense; public int accountId; }
[Serializable] public class CreateCharacterRequest { public string name; public int classId; }
[Serializable] public class ErrorDto { public string message; }
[Serializable] class ClassList { public CharacterClassDto[] items; }
[Serializable] class CharacterList { public CharacterDto[] items; }

public static class ApiClient
{
    public const string BaseUrl = "http://localhost:5099";

    public static IEnumerator Login(string user, string pass, Action<LoginResponse> ok, Action<string> fail)
        => Send(Post("/api/auth/login", JsonUtility.ToJson(new LoginRequest { username = user, password = pass })), null, ok, fail);

    public static IEnumerator GetMe(string token, Action<AccountDto> ok, Action<string> fail)
        => Send(UnityWebRequest.Get(BaseUrl + "/api/accounts/me"), token, ok, fail);

    public static IEnumerator GetClasses(Action<List<CharacterClassDto>> ok, Action<string> fail)
        => SendRaw(UnityWebRequest.Get(BaseUrl + "/api/classes"), null,
            json => ok(new List<CharacterClassDto>(JsonUtility.FromJson<ClassList>("{\"items\":" + json + "}").items)), fail);

    public static IEnumerator GetCharacters(string token, Action<List<CharacterDto>> ok, Action<string> fail)
        => SendRaw(UnityWebRequest.Get(BaseUrl + "/api/characters"), token,
            json => ok(new List<CharacterDto>(JsonUtility.FromJson<CharacterList>("{\"items\":" + json + "}").items)), fail);

    public static IEnumerator CreateCharacter(string token, string name, int classId, Action<CharacterDto> ok, Action<string> fail)
        => Send(Post("/api/characters", JsonUtility.ToJson(new CreateCharacterRequest { name = name, classId = classId })), token, ok, fail);

    public static IEnumerator LevelUp(string token, int id, Action<CharacterDto> ok, Action<string> fail)
        => Send(Post("/api/characters/" + id + "/level-up", ""), token, ok, fail);

    static UnityWebRequest Post(string path, string json)
        => UnityWebRequest.Post(BaseUrl + path, json, "application/json");

    static IEnumerator Send<T>(UnityWebRequest req, string token, Action<T> ok, Action<string> fail)
        => SendRaw(req, token, json => ok(JsonUtility.FromJson<T>(json)), fail);

    static IEnumerator SendRaw(UnityWebRequest req, string token, Action<string> ok, Action<string> fail)
    {
        if (!string.IsNullOrEmpty(token)) req.SetRequestHeader("Authorization", "Bearer " + token);
        req.timeout = 15;

        using (req)
        {
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                ok(req.downloadHandler.text);
                yield break;
            }

            string msg = req.error;
            string body = req.downloadHandler != null ? req.downloadHandler.text : "";
            if (!string.IsNullOrEmpty(body))
            {
                try
                {
                    var err = JsonUtility.FromJson<ErrorDto>(body);
                    if (err != null && !string.IsNullOrEmpty(err.message)) msg = err.message;
                }
                catch (Exception) { /* body không phải JSON lỗi chuẩn */ }
            }
            fail(msg);
        }
    }
}
