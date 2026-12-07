# Pendientes para el Integrante 1

> Resuelto en la integración con la versión del Integrante 1. Los pendientes vigentes están en `PENDIENTES.md`.

## Control del robot en 3D (niveles 3 y 4)

**Estado:** pendiente. Detectado al jugar la build integrada. Archivo: `Assets/Integrante1/Scripts/PlayerController.cs`.

### Qué pasa
El robot cuesta mucho de controlar en 3D y no se pudo probar la caída al vacío.

### Por qué (según el código actual, rama `else` de `FixedUpdate`)
- W/S y A/D aplican torque relativo sin límite de ángulo.
- Al soltar las teclas el robot **no vuelve a la vertical** (en 2.5D sí, con `tiltControl2D`).
- Como los giros son relativos a la inclinación actual, el robot se va torciendo.
- Apoyado en el suelo (`IsGrounded`) las entradas se ponen en cero: no se puede ni girar.

### Propuesta (a decidir por el Integrante 1)
- W/S inclinan hasta un ángulo máximo y el robot se endereza solo al soltar, como en 2.5D.
- A/D giran sobre el eje vertical del mundo, también estando en el suelo.

### Para darlo por resuelto
- Al soltar las teclas el robot queda derecho.
- Se puede girar parado en el suelo.
- Se pueden recorrer los niveles 3 y 4 hasta el portal.
- Al caer al vacío aparece "Sistema caído" y "Reintentar" devuelve vidas y combustible.
- La cámara (`CameraFollow`) sigue el giro sin saltos.
