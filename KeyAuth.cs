using System;
using System.Management;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

public static class KeyAuth
{
    // IMPORTANT: Change this URL to your public server address when you deploy it.
    private static readonly string ApiEndpoint = "http://localhost:3000/verify-key";

    private static string _hwid = null;

    /// <summary>
    /// Gets a unique, stable hardware identifier for the machine.
    /// </summary>
    /// <returns>A unique SHA256 hash representing the machine's hardware.</returns>
    private static string GetHardwareId()
    {
        if (_hwid != null)
        {
            return _hwid;
        }

        try
        {
            // Combine identifiers from CPU and Motherboard for stability
            string cpuId = string.Empty;
            string motherboardId = string.Empty;

            using (var managementObjectSearcher = new ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor"))
            {
                foreach (var mo in managementObjectSearcher.Get())
                {
                    cpuId = mo["ProcessorId"].ToString();
                    break; // Usually only one processor ID
                }
            }

            using (var managementObjectSearcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BaseBoard"))
            {
                foreach (var mo in managementObjectSearcher.Get())
                {
                    motherboardId = mo["SerialNumber"].ToString();
                    break;
                }
            }

            string combinedId = $"{cpuId}-{motherboardId}";

            // Hash the combined string to create a unique, fixed-length identifier
            using (var sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(combinedId));
                _hwid = BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
            }
        }
        catch (Exception ex)
        {
            // Fallback in case WMI fails (e.g., permissions)
            Console.WriteLine($"Error getting HWID: {ex.Message}");
            _hwid = "failed_to_get_hwid";
        }

        return _hwid;
    }

    /// <summary>
    /// Verifies a license key against the remote authentication server.
    /// </summary>
    /// <param name="key">The license key to verify.</param>
    /// <returns>True if the key is valid, false otherwise.</returns>
    public static async Task<bool> VerifyKeyRemotely(string key)
    {
        string hwid = GetHardwareId();

        using (var client = new HttpClient())
        {
            try
            {
                var payload = new { key, hwid };
                var jsonPayload = Newtonsoft.Json.JsonConvert.SerializeObject(payload); // You might need to add the Newtonsoft.Json NuGet package
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json
");

                HttpResponseMessage response = await client.PostAsync(ApiEndpoint, content);
                
                string responseBody = await response.Content.ReadAsStringAsync();
                dynamic result = Newtonsoft.Json.JsonConvert.DeserializeObject(responseBody);

                return result.success;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"API Error: {ex.Message}");
                return false; // Fail safely if the server can't be reached
            }
        }
    }
}

/*
EXAMPLE USAGE IN YOUR APPLICATION:

public async void OnLoginButtonClick(string userEnteredKey)
{
    bool isKeyValid = await KeyAuth.VerifyKeyRemotely(userEnteredKey);

    if (isKeyValid)
    {
        // Unlock the main features of Mellow Aim
        MessageBox.Show("Successfully authenticated!");
        // Proceed to the main application window
    }
    else
    {
        // Show an error message
        MessageBox.Show("Invalid key or key is used on another computer.");
    }
}

*/
