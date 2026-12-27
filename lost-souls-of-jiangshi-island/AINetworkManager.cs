using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

public class PythonClient : MonoBehaviour
{
    private Thread clientThread;
    private TcpClient socketConnection;

    void Start()
    {
        clientThread = new Thread(new ThreadStart(ConnectToPythonServer));
        clientThread.IsBackground = true;
        clientThread.Start();
    }

    private void ConnectToPythonServer()
    {
        try
        {
            socketConnection = new TcpClient("127.0.0.1", 65432);
            Debug.Log("Successfully connected to Python server!");

            SendMessageToServer("Hello from Unity!");

            using (NetworkStream stream = socketConnection.GetStream())
            {
                byte[] buffer = new byte[1024];
                int bytesRead;

                while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) != 0)
                {
                    string incomingMessage = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    Debug.Log("Received from Python server: " + incomingMessage);
                }
            }
        }
        catch (SocketException socketException)
        {
            Debug.LogError("Socket exception: " + socketException);
        }
    }

    public void SendMessageToServer(string message)
    {
        if (socketConnection == null || !socketConnection.Connected)
        {
            Debug.LogWarning("Cannot send message. Not connected to server.");
            return;
        }

        try
        {
            NetworkStream stream = socketConnection.GetStream();
            if (stream.CanWrite)
            {
                byte[] clientMessageAsByteArray = Encoding.UTF8.GetBytes(message);
                stream.Write(clientMessageAsByteArray, 0, clientMessageAsByteArray.Length);
                Debug.Log("Sent to Python server: " + message);
            }
        }
        catch (SocketException socketException)
        {
            Debug.LogError("Socket exception while sending: " + socketException);
        }
    }

    void OnApplicationQuit()
    {
        if (socketConnection != null)
        {
            socketConnection.Close();
        }
        if (clientThread != null && clientThread.IsAlive)
        {
            clientThread.Abort();
        }
    }
}
