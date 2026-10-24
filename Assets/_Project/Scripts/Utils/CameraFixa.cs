using UnityEngine;

/// Camera fixa: olha para o centro da estufa com inclinacao de 'angulo' graus.
/// Coloque na Main Camera (tag MainCamera).
public class CameraFixa : MonoBehaviour
{
    [SerializeField] Vector3 centro = Vector3.zero;
    [SerializeField, Range(10f, 80f)] float angulo = 30f;
    [SerializeField] float distancia = 14f;

    void Start() { Aplicar(); }
    void OnValidate() { Aplicar(); }

    void Aplicar()
    {
        transform.rotation = Quaternion.Euler(angulo, 0f, 0f);
        transform.position = centro - transform.forward * distancia;
    }
}
