using UnityEngine;

public class EnemyMeshChanger : MonoBehaviour
{
    [SerializeField] private GameObject _flyModel;   
    [SerializeField] private GameObject _stayModel;

    private bool defeated;

    private void Awake()
    {
        _flyModel.SetActive(false);
        _stayModel.SetActive(true);
    }
    public void SwitchMesh()
    {
        _stayModel.SetActive(false);
        _flyModel.SetActive(true);
    }
}
