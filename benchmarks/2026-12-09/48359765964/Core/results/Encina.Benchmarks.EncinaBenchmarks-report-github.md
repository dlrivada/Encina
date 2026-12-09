```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.76GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                    | Mean     | Error    | StdDev    | Gen0   | Allocated |
|------------------------------------------ |---------:|---------:|----------:|-------:|----------:|
| Publish_Notification_WithMultipleHandlers | 3.135 μs | 1.593 μs | 0.0873 μs | 0.0458 |   3.75 KB |
| Send_Command_WithInstrumentation          | 3.683 μs | 1.394 μs | 0.0764 μs | 0.0534 |   4.53 KB |
