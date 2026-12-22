```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.278 ns |   5.0470 ns |  0.2766 ns |  0.78 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.546 ns |   0.9066 ns |  0.0497 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.125 ns |   0.0022 ns |  0.0001 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,595.633 ns |  91.5696 ns |  5.0192 ns | 60.95 |    0.40 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    42.587 ns |   5.6316 ns |  0.3087 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,947.311 ns | 317.9543 ns | 17.4281 ns | 45.73 |    0.46 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,702.190 ns |  32.8213 ns |  1.7990 ns | 63.45 |    0.40 | 0.1564 |    2680 B |          NA |
