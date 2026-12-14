using System.Linq;
using NUnit.Framework;
using Unit404.Integrante4.Core;

// Requisito 8 del curso (GDD 13): los creditos muestran los nombres completos de los cuatro integrantes.
public class CreditosTests
{
    static readonly string[] Integrantes =
    {
        "Edysson Darwin Quispe Marca",
        "Victor Gonzalo Maldonado Vilca",
        "Benjamin Mamani Cespedes",
        "Victor Narciso Mamani Anahua",
    };

    [Test]
    public void LosCreditos_TienenLosNombresCompletosDelEquipo()
    {
        string todo = string.Join("\n", StoryScripts.Credits);
        foreach (string n in Integrantes)
            Assert.IsTrue(todo.Contains(n), "falta en los creditos: " + n);
    }

    [Test]
    public void CadaNombre_VaEnSuPropiaLinea()
    {
        foreach (string n in Integrantes)
            Assert.AreEqual(1, StoryScripts.Credits.Count(l => l.Contains(n)), n);
    }
}
