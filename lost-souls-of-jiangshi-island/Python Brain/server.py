import socket

HOST = '127.0.0.1'  
PORT = 65432        

server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)

server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)

server.bind((HOST, PORT))
server.listen(1)
print(f"Python Server is up! Waiting for Unity on port {PORT}...")

try:
    client_socket, client_address = server.accept()
    print(f"Unity successfully connected from: {client_address}")

    while True:
        data = client_socket.recv(1024)
        if not data:
            print("Unity closed the connection.")
            break
            
        print(f"Received from Unity: {data.decode('utf-8')}")
        
except KeyboardInterrupt:
    print("\nShutting down server manually.")
finally:
    server.close()
