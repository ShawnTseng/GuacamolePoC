# GuacamolePoC

A proof-of-concept .NET application demonstrating direct integration with Apache Guacamole's `guacd` daemon for remote desktop protocol (RDP) connections.

## 📋 Overview

This project showcases how to programmatically connect to Apache Guacamole's proxy daemon (`guacd`) using C#, bypassing the traditional web interface. It implements the Guacamole protocol handshake and establishes RDP connections to remote servers.

## 🎯 Features

- **Direct guacd Integration**: Communicates directly with guacd daemon via TCP socket (port 4822)
- **RDP Connection Support**: Establishes secure RDP connections with NLA authentication
- **Protocol Handshake Implementation**: Implements the complete Guacamole protocol handshake sequence
- **Docker Compose Setup**: Includes ready-to-use Docker configuration for guacd and Guacamole web interface
- **Custom Protocol Client**: Parses and generates Guacamole protocol instructions

## 🏗️ Architecture

```
┌─────────────────┐       TCP:4822        ┌──────────┐      RDP:3391      ┌─────────────┐
│  .NET Console   │ ──────────────────►   │  guacd   │ ──────────────────►│ RDP Server  │
│  Application    │  Guacamole Protocol   │  Daemon  │  Remote Desktop    │ (Azure VM)  │
└─────────────────┘                       └──────────┘                    └─────────────┘
```

## 📁 Project Structure

```
GuacamolePoC/
├── Program.cs                 # Main entry point with handshake logic
├── GuacamoleProxyClient.cs   # TCP client for guacd communication
├── docker-compose.yml        # Docker setup for guacd + web UI
├── user-mapping.xml          # Guacamole web UI user configuration
├── GuacamolePoC.csproj       # .NET 10.0 project file
└── README.md                 # This file
```

## 🚀 Getting Started

### Prerequisites

- **.NET SDK 10.0** or later
- **Docker** and **Docker Compose**
- **Remote RDP Server** (Windows Server or Desktop with RDP enabled)

### Installation

1. **Clone or navigate to the project directory**:
   ```bash
   cd d:\_playground\GuacamolePoC
   ```

2. **Start the Guacamole services** using Docker Compose:
   ```bash
   docker-compose up -d
   ```

   This will start:
   - `guacd` on port 4822 (proxy daemon)
   - `guacamole-web` on port 8080 (web interface)

3. **Verify services are running**:
   ```bash
   docker ps
   ```

### Configuration

Edit the connection parameters in [Program.cs](Program.cs):

```csharp
var config = new Dictionary<string, string>
{
    { "hostname", "YOUR_SERVER_IP" },    // Target RDP server
    { "port", "3389" },                  // RDP port (default: 3389)
    { "username", "YOUR_USERNAME" },     // RDP username
    { "password", "YOUR_PASSWORD" },     // RDP password
    { "ignore-cert", "true" },           // Ignore certificate warnings
    { "security", "nla" },               // Security mode (nla/tls/any)
    { "width", "1024" },                 // Screen width
    { "height", "768" },                 // Screen height
    { "dpi", "96" }                      // DPI setting
};
```

### Running the Application

```bash
dotnet run
```

**Expected output**:
```
[*] Connecting to guacd at 127.0.0.1:4822...
[*] Connected to guacd.
-> Sent: 6.select,3.rdp;
<- Recv: 4.args,8.hostname,4.port,...;
-> Sent: 4.size,4.1024,3.768,2.96;
-> Sent: 7.connect,12.20.59.13.107,4.3391,...;
<- Recv: 5.ready,36.xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx;
✅ Handshake Successful! Connection ID: xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx
```

## 🔧 How It Works

### Guacamole Protocol Handshake

The application implements the 4-step handshake sequence:

1. **Select Protocol**: Client sends `select,rdp;`
2. **Receive Args**: guacd responds with supported parameter list
3. **Send Connect**: Client sends connection parameters in correct order
4. **Receive Ready**: guacd confirms connection with unique ID

### Protocol Format

Guacamole protocol uses length-prefixed strings:

```
<length>.<value>,<length>.<value>,...;
```

Example:
```
6.select,3.rdp;
```

## 🌐 Accessing Web Interface

While the console app demonstrates programmatic access, you can also use the web interface:

1. **Navigate to**: http://localhost:8080/guacamole
2. **Login credentials**:
   - Username: `admin`
   - Password: `password`
3. **Select**: "Test RDP Server" connection

## 📚 Key Components

### GuacamoleProxyClient

A custom TCP client that:
- Connects to guacd daemon
- Encodes/decodes Guacamole protocol instructions
- Handles async socket communication

**Key Methods**:
- `ConnectAsync()`: Establishes TCP connection
- `SendInstructionAsync()`: Sends formatted protocol instructions
- `ReadInstructionAsync()`: Reads and parses protocol responses

### Program.cs

Implements the connection workflow:
- Configures RDP connection parameters
- Executes handshake sequence
- Parses parameter arguments
- Validates connection success

## 🛠️ Customization

### Adding New Parameters

Extend the `config` dictionary in [Program.cs](Program.cs):

```csharp
{ "color-depth", "32" },
{ "enable-audio", "true" },
{ "enable-printing", "true" }
```

### Supporting Other Protocols

Change the protocol in the select instruction:

```csharp
await proxy.SendInstructionAsync("select", "vnc");  // VNC
await proxy.SendInstructionAsync("select", "ssh");  // SSH
await proxy.SendInstructionAsync("select", "rdp");  // RDP
```

## 📦 Docker Services

### guacd (Proxy Daemon)
- **Image**: `guacamole/guacd:1.5.4`
- **Port**: 4822
- **Purpose**: Handles protocol translation and remote connections

### guacamole-web (Web Interface)
- **Image**: `guacamole/guacamole:1.5.4`
- **Port**: 8080
- **Purpose**: Provides browser-based remote desktop access

## 🔍 Troubleshooting

### Connection Refused
```
docker ps
```
Ensure guacd container is running on port 4822

### Authentication Failed
- Verify RDP credentials in config
- Check `security` parameter matches server requirements
- Try setting `security` to `"any"` for testing

### Certificate Errors
- Set `"ignore-cert"` to `"true"` for self-signed certificates
- For production, properly configure SSL certificates

### Port Conflicts
If port 4822 or 8080 is in use, modify [docker-compose.yml](docker-compose.yml):
```yaml
ports:
  - "14822:4822"  # Change host port
```

## 🔐 Security Considerations

⚠️ **This is a proof-of-concept**. For production use:

- Remove hardcoded credentials from source code
- Use environment variables or secure configuration
- Implement proper authentication/authorization
- Enable SSL/TLS for guacd connections
- Validate and sanitize all user inputs
- Use secure credential storage (Azure Key Vault, etc.)

## 📖 References

- [Apache Guacamole Documentation](https://guacamole.apache.org/doc/gug/)
- [Guacamole Protocol Reference](https://guacamole.apache.org/doc/gug/protocol.html)
- [guacd Documentation](https://guacamole.apache.org/doc/gug/guacamole-architecture.html#guacd)

## 🧪 Testing

To test the web interface connection independently:
```bash
# Access web UI
http://localhost:8080/guacamole

# Login: admin / password
# Connect to "Test RDP Server"
```

## 📝 License

This is a proof-of-concept project for educational purposes.

## 👥 Contributing

This is a PoC project. Feel free to fork and extend for your use cases.

## 🏷️ Version

- **.NET**: 10.0
- **Guacamole**: 1.5.4
- **Docker Compose**: v3

---

**Note**: Remember to update the RDP server credentials in both [Program.cs](Program.cs) and [user-mapping.xml](user-mapping.xml) before running.
