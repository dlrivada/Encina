```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.5692 ns |    19.6284 ns |  1.0759 ns |  0.89 |    0.04 |      - |         - |          NA |
| TypeCheck_Cached               |    11.3524 ns |     2.1172 ns |  0.1160 ns |  0.30 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9393 ns |     0.1670 ns |  0.0092 ns |  0.02 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,916.5427 ns |   118.2226 ns |  6.4802 ns | 50.65 |    1.95 | 0.0305 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    37.8869 ns |    31.4182 ns |  1.7221 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,567.4889 ns | 1,117.4906 ns | 61.2534 ns | 41.43 |    2.12 | 0.0229 |    2064 B |          NA |
| Send_Query_CacheHit            | 1,999.5257 ns |   259.3118 ns | 14.2138 ns | 52.85 |    2.05 | 0.0305 |    2680 B |          NA |
