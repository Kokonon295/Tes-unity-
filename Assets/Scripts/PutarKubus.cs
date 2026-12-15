using UnityEngine;

// Script tes: kubus berputar + teks di layar, bukti APK Unity jalan di HP.
public class PutarKubus : MonoBehaviour
{
    private void Update()
    {
        transform.Rotate(0f, 60f * Time.deltaTime, 30f * Time.deltaTime);
        float s = 1f + 0.15f * Mathf.Sin(Time.time * 2f);
        transform.localScale = new Vector3(s, s, s);
    }

    private void OnGUI()
    {
        GUI.skin.label.fontSize = 56;
        GUI.skin.label.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(0, 40, Screen.width, 120), "Tes Unity jalan!");
    }
}
