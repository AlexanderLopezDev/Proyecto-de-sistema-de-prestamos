using MySqlConnector;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace Aplicacion_De_Prestamo
{
    public partial class frmLogin : Form
    {
        public frmLogin()
        {
            InitializeComponent();
        }

        private void lnkTogglePassword_LinkClicked(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
            lnkTogglePassword.Text = txtPassword.UseSystemPasswordChar ? "Mostrar" : "Ocultar";
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            String usuario = txtUsuario.Text.Trim();
            String contraseña = txtPassword.Text;

            if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(contraseña))
            {
                MessageBox.Show("Por favor, ingrese usuario y contraseña", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string connectionString = "Server=localhost;Database=prestamos_db;User ID=root;Password=Jando0912/;";

            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();

                    string query = "SELECT rol FROM usuarios WHERE nombre = @nombre AND contrasena = @contrasena";

                    using (var command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@nombre", usuario);
                        command.Parameters.AddWithValue("@contrasena", contraseña);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string rol = reader.GetString("rol");

                                if (rol == "admin")
                                {
                                    MessageBox.Show("Bienvenido, tienes acceso de administrador", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                }
                                else 
                                {
                                    MessageBox.Show("Bienvenido, tienes acceso de usuario", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                }
                            }
                            else
                            {
                                MessageBox.Show("Usuario o contraseña incorrectos", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                }
            }
                catch (MySqlException ex)
            {
                MessageBox.Show("Error al conectar a la base de datos: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }
    }
}
