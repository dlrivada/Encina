```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    32.212 ns |   1.8477 ns |  0.1013 ns |  0.82 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    12.075 ns |   0.3576 ns |  0.0196 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.005 ns |   0.0890 ns |  0.0049 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,038.760 ns |  66.3984 ns |  3.6395 ns | 51.95 |    0.09 | 0.0305 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    39.246 ns |   0.7022 ns |  0.0385 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,591.629 ns |  89.1854 ns |  4.8886 ns | 40.56 |    0.11 | 0.0229 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,089.865 ns | 189.3016 ns | 10.3763 ns | 53.25 |    0.23 | 0.0305 |    2680 B |          NA |
