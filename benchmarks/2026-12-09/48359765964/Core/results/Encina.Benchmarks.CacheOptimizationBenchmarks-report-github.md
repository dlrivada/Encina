```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    46.317 ns |   6.2467 ns |  0.3424 ns |  0.94 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.014 ns |   0.5641 ns |  0.0309 ns |  0.30 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.308 ns |   0.1563 ns |  0.0086 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,623.260 ns | 206.1792 ns | 11.3014 ns | 73.34 |    0.60 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    49.404 ns |   8.0694 ns |  0.4423 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,723.485 ns | 208.9177 ns | 11.4515 ns | 55.13 |    0.47 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,658.339 ns | 313.2469 ns | 17.1701 ns | 74.05 |    0.65 | 0.1564 |    2680 B |          NA |
