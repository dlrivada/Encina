```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    42.088 ns |  14.1805 ns |  0.7773 ns |  0.84 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.330 ns |   0.2404 ns |  0.0132 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.303 ns |   0.0240 ns |  0.0013 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,538.506 ns | 150.4004 ns |  8.2440 ns | 70.59 |    0.39 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    50.125 ns |   5.3603 ns |  0.2938 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,782.562 ns | 161.0772 ns |  8.8292 ns | 55.51 |    0.32 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,697.730 ns | 539.2870 ns | 29.5601 ns | 73.77 |    0.63 | 0.1564 |    2680 B |          NA |
