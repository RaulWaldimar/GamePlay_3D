using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class CinematicaVideo : MonoBehaviour
{
    [Header("Escena siguiente")]
    public string siguienteEscena = "Escena1";

    [Header("Opciones")]
    public bool permitirSaltar = true;
    public float tiempoEsperaSinVideo = 1.5f;

    private VideoPlayer videoPlayer;
    private bool cargandoSiguiente;

    void Start()
    {
        videoPlayer = GetComponent<VideoPlayer>();

        // Aplicar volumen global configurado desde Menu_inicio
        float volumen = PlayerPrefs.GetFloat("MasterVolume", AudioListener.volume);
        AudioListener.volume = Mathf.Clamp01(volumen);

        if (videoPlayer == null)
        {
            CargarSiguienteEscena();
            return;
        }

        if (videoPlayer.audioOutputMode == VideoAudioOutputMode.Direct)
        {
            for (ushort i = 0; i < videoPlayer.controlledAudioTrackCount; i++)
                videoPlayer.SetDirectAudioVolume(i, AudioListener.volume);
        }

        videoPlayer.loopPointReached += AlTerminarVideo;
        videoPlayer.errorReceived += AlOcurrirErrorVideo;

        if (videoPlayer.clip == null && string.IsNullOrEmpty(videoPlayer.url))
        {
            Debug.LogWarning("[CinematicaVideo] No hay VideoClip válido asignado. Avanzando a " + siguienteEscena);
            Invoke(nameof(CargarSiguienteEscena), tiempoEsperaSinVideo);
            return;
        }

        if (!videoPlayer.isPlaying)
            videoPlayer.Play();
    }

    void Update()
    {
        if (cargandoSiguiente || !permitirSaltar) return;

        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.Escape))
        {
            CargarSiguienteEscena();
        }
    }

    void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= AlTerminarVideo;
            videoPlayer.errorReceived -= AlOcurrirErrorVideo;
        }
    }

    private void AlTerminarVideo(VideoPlayer vp)
    {
        CargarSiguienteEscena();
    }

    private void AlOcurrirErrorVideo(VideoPlayer vp, string message)
    {
        Debug.LogWarning("[CinematicaVideo] Error al reproducir video: " + message + ". Avanzando a " + siguienteEscena);
        CargarSiguienteEscena();
    }

    public void CargarSiguienteEscena()
    {
        if (cargandoSiguiente) return;
        cargandoSiguiente = true;
        SceneManager.LoadScene(siguienteEscena);
    }
}
