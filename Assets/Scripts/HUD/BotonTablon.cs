using UnityEngine;
using UnityEngine.EventSystems;

// Brillo dorado y un poco más grande al pasar el ratón o seleccionar con teclado.
public class BotonTablon : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public GameObject brillo;
    public float escalaEncima = 1.04f;

    Vector3 escalaBase = Vector3.one;

    void Awake() => escalaBase = transform.localScale;
    void OnEnable() => Marcar(false);
    public void OnPointerEnter(PointerEventData e) => Marcar(true);
    public void OnPointerExit(PointerEventData e) => Marcar(false);
    public void OnSelect(BaseEventData e) => Marcar(true);
    public void OnDeselect(BaseEventData e) => Marcar(false);

    void Marcar(bool encima)
    {
        if (brillo) brillo.SetActive(encima);
        transform.localScale = escalaBase * (encima ? escalaEncima : 1f);
    }
}
