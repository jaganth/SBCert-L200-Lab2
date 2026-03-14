using Azure.Identity;
using Azure.Messaging.ServiceBus;
using System;
using System.Threading.Tasks;

namespace SendReceiveQueue
{
    class Program
    {
        // Configuration - Service Bus namespace URL (without connection string)
        // Format: https://<your-namespace>.servicebus.windows.net or sb://<your-namespace>.servicebus.windows.net
        static string fullyQualifiedNamespace = "[REPLACE-WITH-NAMESPACE-URL]"; // e.g., "myservicebus.servicebus.windows.net"
        static string queueName = "SBLab2Queue";

        static void Main(string[] args)
        {
            MainAsync().GetAwaiter().GetResult();
        }

        static async Task MainAsync()
        {
            try
            {
                // Create a ServiceBusClient that uses Managed Identity (DefaultAzureCredential)
                // DefaultAzureCredential will automatically use the appropriate credentials:
                // - Managed Identity if running in Azure (App Service, Function App, Container Apps, etc.)
                // - Azure CLI credentials if you're authenticated locally
                // - Environment variables if set
                // - Interactive login as a fallback
                var client = new ServiceBusClient(fullyQualifiedNamespace, new DefaultAzureCredential());

                // Create a sender to send messages to the queue
                var sender = client.CreateSender(queueName);

                // Create a receiver and processor to handle messages
                var processor = client.CreateProcessor(queueName, new ServiceBusProcessorOptions
                {
                    AutoCompleteMessages = false,
                    MaxConcurrentCalls = 1
                });

                // Set up the message handler
                processor.ProcessMessageAsync += ProcessMessageHandler;
                processor.ProcessErrorAsync += ProcessErrorHandler;

                // Start processing messages
                await processor.StartProcessingAsync();

                // Send 3 messages to the queue
                Console.WriteLine("Sending Message 1");
                await sender.SendMessageAsync(new ServiceBusMessage("Hello World!") { MessageId = "deadbeef-dead-beef-dead-beef00000075" });
                Console.WriteLine("Sending Message 2");
                await sender.SendMessageAsync(new ServiceBusMessage("Hello World!") { MessageId = "deadbeef-dead-beef-dead-beef00000075" });
                Console.WriteLine("Sending Message 3");
                await sender.SendMessageAsync(new ServiceBusMessage("Hello World!") { MessageId = "deadbeef-dead-beef-dead-beef00000075" });

                // Wait for keypress or timeout (30 seconds)
                await Task.WhenAny(
                    Task.Run(() => Console.ReadKey()),
                    Task.Delay(TimeSpan.FromSeconds(30))
                );

                // Stop processing
                await processor.StopProcessingAsync();

                // Clean up resources
                await sender.DisposeAsync();
                await processor.DisposeAsync();
                await client.DisposeAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine($"Details: {ex}");
            }
        }

        // Handler to process messages
        static async Task ProcessMessageHandler(ProcessMessageEventArgs args)
        {
            try
            {
                // Trace out the MessageId property of received message
                Console.WriteLine($"Receiving message - {args.Message.MessageId}");

                // Complete the message - remove it from the queue
                await args.CompleteMessageAsync(args.Message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing message: {ex.Message}");
                // Abandon the message to return it to the queue
                await args.AbandonMessageAsync(args.Message);
            }
        }

        // Handler for processing errors
        static async Task ProcessErrorHandler(ProcessErrorEventArgs args)
        {
            Console.WriteLine($"Error: {args.Exception.Message}");
            await Task.CompletedTask;
        }
    }
}
