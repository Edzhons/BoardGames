using UnityEngine;
using System.Collections;

public class SetActiveScript : MonoBehaviour

{
    public GameObject window2;

    public void ToggleActiveAfterDelay(float delay)

    {
        if (!gameObject.activeInHierarchy)
        {
            if (window2 != null)
                window2.SetActive(false);
            gameObject.SetActive(true);
            return;
        }

        StartCoroutine(ToggleActiveCoroutine(delay));
    }

    private IEnumerator ToggleActiveCoroutine(float delay)

    {
        yield return new WaitForSeconds(delay);
        window2.SetActive(!window2.activeSelf);
        gameObject.SetActive(!gameObject.activeSelf);
    }

}
