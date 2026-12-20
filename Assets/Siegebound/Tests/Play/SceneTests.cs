using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;
using System.Collections;
public class SceneTests
{
    [UnityTest]
    public IEnumerator BattlefieldStarts()
    {
        yield return SceneManager.LoadSceneAsync("Battlefield");
        yield return null;
        yield return null;
        Assert.IsNotNull(GameObject.Find("Battlefield").GetComponent<Camera>());
        Assert.IsTrue(Resources.Load<Shader>("Diorama").isSupported);
    }
}
