using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class ConnectUiScript : MonoBehaviour
{
    [SerializeField] private Button hostbutton;
    [SerializeField] private Button clientbutton;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        hostbutton.onClick.AddListener(HostButtonOnClick);
        clientbutton.onClick.AddListener(ClientButtonOnClick);
    }

    private void HostButtonOnClick()
    {
        NetworkManager.Singleton.StartHost();
    }

    private void ClientButtonOnClick()
    {
        NetworkManager.Singleton.StartClient();
    }
}
