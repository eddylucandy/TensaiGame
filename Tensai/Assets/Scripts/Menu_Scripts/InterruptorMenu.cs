using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Toggle))]
public sealed class InterruptorMenu : MonoBehaviour
{
    [SerializeField] RectTransform interruptor;

    void OnEnable()
    {
        Toggle control = GetComponent<Toggle>();
        control.onValueChanged.AddListener(Mostrar);
        Mostrar(control.isOn);
    }

    void OnDisable() => GetComponent<Toggle>().onValueChanged.RemoveListener(Mostrar);

    void Mostrar(bool activo)
    {
        if (interruptor) interruptor.localScale = new Vector3(activo ? 1 : -1, 1, 1);
    }
}
