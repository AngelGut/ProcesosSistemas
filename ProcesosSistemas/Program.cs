// ------------------------------------------------------------
// Simulador básico de SO: Productor-Consumidor (Consola C#)
// - Cola compartida con capacidad fija (buffer)
// - Semáforos para contar espacios vacíos/llenos
// - lock para exclusión mutua al acceder al buffer
//
// NOTA: Todo el código está explicado en comentarios.
// ------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Threading;

class Program
{
    // ------------------ VARIABLES GLOBALES ------------------

    // Cola que actúa como almacén temporal (buffer compartido)
    static readonly Queue<int> buffer = new Queue<int>();

    // Capacidad máxima del buffer
    static readonly int bufferSize = 5;

    // Semáforo que cuenta "espacios vacíos" disponibles en el buffer
    // Comienza en 'bufferSize' porque inicialmente todo está vacío.
    static readonly SemaphoreSlim empty = new SemaphoreSlim(initialCount: 5);

    // Semáforo que cuenta "elementos disponibles" para consumir
    // Comienza en 0 porque al inicio no hay nada producido.
    static readonly SemaphoreSlim full = new SemaphoreSlim(initialCount: 0);

    // Objeto para exclusión mutua (sección crítica sobre la cola)
    static readonly object lockObject = new object();

    // Cantidad de ítems a producir/consumir (para cerrar la demo)
    static readonly int totalItems = 10;

    // Generador de aleatorios por hilo (evita conflictos con Random compartido)
    static readonly ThreadLocal<Random> rng =
        new ThreadLocal<Random>(() => new Random(unchecked(Environment.TickCount * 31 + Thread.CurrentThread.ManagedThreadId)));

    // ------------------ PUNTO DE ENTRADA ------------------
    static void Main()
    {
        Console.Title = "Simulador de Sistemas Operativos";
        MostrarMenuPrincipal();
    }

    // ------------------ MENÚ PRINCIPAL ------------------
    static void MostrarMenuPrincipal()
    {
        while (true) // bucle para no salir hasta que el usuario lo decida
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("==========================================");
            Console.WriteLine("     SIMULADOR DE SISTEMAS OPERATIVOS");
            Console.WriteLine("==========================================");
            Console.ResetColor();

            Console.WriteLine("Seleccione una opción:\n");
            Console.WriteLine("1. Process Synchronization");
            Console.WriteLine("0. Salir");
            Console.Write("\nOpción: ");

            string? opcion = Console.ReadLine();

            if (opcion == "1")
            {
                MostrarMenuSincronizacion();
            }
            else if (opcion == "0")
            {
                Console.WriteLine("\nSaliendo del simulador...");
                return; // salir del programa
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\nOpción inválida. Presione una tecla para continuar...");
                Console.ResetColor();
                Console.ReadKey(true);
            }
        }
    }

    // ------------------ MENÚ DE SINCRONIZACIÓN ------------------
    static void MostrarMenuSincronizacion()
    {
        while (true)
        {
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("--- Process Synchronization ---\n");
            Console.ResetColor();

            Console.WriteLine("Seleccione un problema:\n");
            Console.WriteLine("1. Productor - Consumidor");
            Console.WriteLine("0. Volver");
            Console.Write("\nOpción: ");

            string? opcion = Console.ReadLine();

            if (opcion == "1")
            {
                EjecutarProductorConsumidor();
            }
            else if (opcion == "0")
            {
                // Volver al menú principal
                return;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\nOpción inválida. Presione una tecla para continuar...");
                Console.ResetColor();
                Console.ReadKey(true);
            }
        }
    }

    // ------------------ EJECUTAR PRODUCTOR-CONSUMIDOR ------------------
    static void EjecutarProductorConsumidor()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("Iniciando simulación: Productor - Consumidor\n");
        Console.ResetColor();

        // Limpiar estado por si el usuario ejecuta varias veces la demo
        lock (lockObject)
        {
            buffer.Clear();
            // reajustar semáforos a su estado inicial
            // (como no hay método "Reset", ajustamos consumiendo/liberando hasta el valor deseado)
        }
        // Aseguramos que 'empty' quede en bufferSize y 'full' en 0
        // (Bloque utilitario)
        SetSemaphoreCount(empty, bufferSize);
        SetSemaphoreCount(full, 0);

        // Crear hilos
        Thread productor = new Thread(Productor) { Name = "Productor" };
        Thread consumidor = new Thread(Consumidor) { Name = "Consumidor" };

        // Arrancar hilos
        productor.Start();
        consumidor.Start();

        // Esperar a que terminen
        productor.Join();
        consumidor.Join();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("\nSimulación terminada correctamente.");
        Console.ResetColor();

        Console.WriteLine("\nPresione una tecla para volver al menú...");
        Console.ReadKey(true);
    }

    // Utilidad para fijar el "conteo" de un SemaphoreSlim a un valor dado
    // Consumimos o liberamos hasta alcanzar 'target'
    static void SetSemaphoreCount(SemaphoreSlim sem, int target)
    {
        // Intentamos aproximarnos soltando permisos si hace falta
        while (sem.CurrentCount < target) sem.Release();
        // O consumiendo si hay de más
        while (sem.CurrentCount > target) sem.Wait(0);
    }

    // ------------------ MÉTODO PRODUCTOR ------------------
    static void Productor()
    {
        for (int i = 1; i <= totalItems; i++)
        {
            int item = rng.Value!.Next(100); // número aleatorio 0..99

            // Espera un espacio libre en el buffer
            empty.Wait();

            // Sección crítica: encolar el item
            lock (lockObject)
            {
                buffer.Enqueue(item);
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[Productor] Produjo: {item} | Buffer: {buffer.Count}/{bufferSize}");
                Console.ResetColor();
            }

            // Indicar que hay un elemento más disponible para consumir
            full.Release();

            // Simular trabajo del productor
            Thread.Sleep(500);
        }
    }

    // ------------------ MÉTODO CONSUMIDOR ------------------
    static void Consumidor()
    {
        for (int i = 1; i <= totalItems; i++)
        {
            // Esperar a que exista al menos un elemento en el buffer
            full.Wait();

            int item;
            // Sección crítica: desencolar el item
            lock (lockObject)
            {
                item = buffer.Dequeue();
                Console.ForegroundColor = ConsoleColor.Magenta;
                Console.WriteLine($"\t[Consumidor] Consumió: {item} | Buffer: {buffer.Count}/{bufferSize}");
                Console.ResetColor();
            }

            // Señalar que quedó un espacio vacío disponible en el buffer
            empty.Release();

            // Simular trabajo del consumidor
            Thread.Sleep(800);
        }
    }
}
