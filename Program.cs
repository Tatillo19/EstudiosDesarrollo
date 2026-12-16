using System;
using System.Collections.Generic;
using System.IO;
using MySql.Data.MySqlClient;

class Program {
    static void Main(string[] args) {
        string rutaCsv = "Data/indie-games-developers.csv";
        string connectionString = "Server=localhost;Database=ESTUDIOSDESARROLLO;User ID=root;Password=admin;";

        // Comprobamos que el archivo exista antes de empezar
        if (!File.Exists(rutaCsv)) {
            Console.WriteLine("No se encuentra el archivo CSV en: " + rutaCsv);
            return;
        }

        string[] lineas = File.ReadAllLines(rutaCsv);
        MySqlConnection connection = new MySqlConnection(connectionString);

        try {
            connection.Open();
            Console.WriteLine("Conectado a MySQL. Importando datos...");

            // Empezamos en 1 para saltar la primera fila de títulos
            for (int i = 1; i < lineas.Length; i++) {
                // Si la línea está vacía, pasamos a la siguiente
                if (lineas[i].Trim() == "") {
                    continue;
                }

                List<string> campos = TrocearLineaCsv(lineas[i]);

                // Cogemos solo los datos que nos interesan (saltamos Area y Notes)
                if (campos.Count >= 5) {
                    string nombreEstudio = campos[0];
                    string ciudad = campos[1];
                    string pais = campos[3];
                    string juegosTexto = campos[4];

                    // 1. Guardamos el estudio en su tabla
                    string queryEstudio = "INSERT INTO ESTUDIO (nombre, ciudad, pais) VALUES (@Nombre, @Ciudad, @Pais)";
                    MySqlCommand cmdEstudio = new MySqlCommand(queryEstudio, connection);
                    cmdEstudio.Parameters.AddWithValue("@Nombre", nombreEstudio);
                    cmdEstudio.Parameters.AddWithValue("@Ciudad", ciudad);
                    cmdEstudio.Parameters.AddWithValue("@Pais", pais);
                    cmdEstudio.ExecuteNonQuery();

                    // Cogemos el ID que MySQL le acaba de dar a este estudio
                    long idEstudio = cmdEstudio.LastInsertedId;

                    // 2. Si tiene juegos, los separamos por comas y los guardamos uno a uno
                    if (juegosTexto != "") {
                        string[] listaJuegos = juegosTexto.Split(',');

                        foreach (string juego in listaJuegos) {
                            string nombreJuego = juego.Trim();
                            if (nombreJuego != "") {
                                string queryJuego = "INSERT INTO VIDEOJUEGO (nombre, id_estudio) VALUES (@Nombre, @IdEstudio)";
                                MySqlCommand cmdJuego = new MySqlCommand(queryJuego, connection);
                                cmdJuego.Parameters.AddWithValue("@Nombre", nombreJuego);
                                cmdJuego.Parameters.AddWithValue("@IdEstudio", idEstudio);
                                cmdJuego.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }

            Console.WriteLine("Importación completada.");
        }
        catch (Exception ex) {
            Console.WriteLine("Error: " + ex.Message);
        }
        finally {
            // Cerramos siempre la conexión al terminar
            connection.Close();
        }
    }

    // Separa los datos por comas sin cortar lo que va entre comillas
    static List<string> TrocearLineaCsv(string linea) {
        List<string> campos = new List<string>();
        string campoActual = "";
        bool dentroDeComillas = false;

        for (int i = 0; i < linea.Length; i++) {
            char c = linea[i];

            if (c == '"') {
                dentroDeComillas = !dentroDeComillas;
            }
            else if (c == ',' && !dentroDeComillas) {
                campos.Add(campoActual.Trim());
                campoActual = "";
            }
            else {
                campoActual += c;
            }
        }

        campos.Add(campoActual.Trim());
        return campos;
    }
}