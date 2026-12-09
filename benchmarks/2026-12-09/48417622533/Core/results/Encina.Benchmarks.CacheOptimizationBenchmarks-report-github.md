```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    45.629 ns |   1.6402 ns |  0.0899 ns |  0.93 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.002 ns |   0.3045 ns |  0.0167 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.307 ns |   0.0921 ns |  0.0050 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,532.086 ns | 207.5551 ns | 11.3768 ns | 71.65 |    0.80 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    49.299 ns |  11.2847 ns |  0.6186 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,533.281 ns | 101.7047 ns |  5.5748 ns | 51.39 |    0.56 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,588.511 ns | 434.6016 ns | 23.8220 ns | 72.80 |    0.89 | 0.1564 |    2680 B |          NA |
