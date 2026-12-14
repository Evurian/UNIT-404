using System.Collections;
using UnityEngine;
using Jefe58 = Unit404.Integrante3.Jefes.JefeBase;

// Sonidos y musica de un jefe 5-8 (lo pone SonidosJefes58): suena cada accion que avisa su JefeBase y
// lleva su musica de tres fases mientras pelea.
public class AudioJefe58 : MonoBehaviour
{
    Jefe58 jefe;
    string nombre;
    MusicaJefe musica;
    float ultimoDano = -10f;

    public string Nombre => nombre;
    public MusicaJefe Musica => musica;
    public string UltimoSonido { get; private set; } = "";

    void Awake()
    {
        jefe = GetComponent<Jefe58>();
        nombre = SonidosJefes58.Nombre(jefe);
        if (nombre.Length == 0) return;
        musica = MusicaJefe.Crear(jefe, nombre, SonidosI2.Clip(nombre + "_musica"), SonidosI2.Clip(nombre + "_musica_fase2"),
            SonidosI2.Clip(nombre + "_musica_fase3"), SonidosJefes58.VolumenMusica);
    }

    void Update()
    {
        if (musica == null || jefe == null) return;
        musica.Fase(jefe.Fase);
        musica.Sonar(jefe.Activo && !jefe.Derrotado);
    }

    public void Accion(string accion, Vector3 donde, float espera)
    {
        if (nombre.Length == 0) return;
        string clave = SonidosJefes58.Clave(accion);
        if (clave == "dano" || clave == "dano_directo")
        {
            if (clave == "dano" && Time.time - ultimoDano < SonidosJefes58.SeparacionDano) return;
            ultimoDano = Time.time;
        }
        if (clave == "peligro")
        {
            Sonar("peligro_aviso", donde);
            if (isActiveAndEnabled) StartCoroutine(Despues(Mathf.Max(0f, espera), "peligro_golpe", donde));
            return;
        }
        Sonar(clave, donde);
    }

    void Sonar(string clave, Vector3 donde)
    {
        AudioClip c = SonidosI2.Clip(nombre + "_" + clave);
        if (c == null) return;
        UltimoSonido = c.name;
        SonidosI2.Reproducir(c, donde);
    }

    IEnumerator Despues(float s, string clave, Vector3 donde)
    {
        yield return new WaitForSeconds(s);
        Sonar(clave, donde);
    }
}
