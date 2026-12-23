using UnityEngine;
using UnityEngine.SceneManagement;

public class BattleStarter : MonoBehaviour {
    [SerializeField]
    BatallionSO allies;

    [SerializeField]
    BatallionSO enemies;

    void Start() {
        BattleSession.Set(allies, enemies);
        SceneManager.LoadScene("Battle");
    }
}
