```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    32.244 ns |   0.2751 ns | 0.0151 ns |  0.82 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    11.988 ns |   0.2909 ns | 0.0159 ns |  0.31 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.006 ns |   0.0685 ns | 0.0038 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,030.901 ns | 142.7984 ns | 7.8273 ns | 51.74 |    0.34 | 0.0305 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    39.254 ns |   4.6675 ns | 0.2558 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,513.516 ns |  75.9322 ns | 4.1621 ns | 38.56 |    0.24 | 0.0229 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,054.117 ns |  87.9380 ns | 4.8202 ns | 52.33 |    0.31 | 0.0305 |    2680 B |          NA |
