```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    34.230 ns |     5.1849 ns |  0.2842 ns |  0.80 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    11.692 ns |     2.7450 ns |  0.1505 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.125 ns |     0.0044 ns |  0.0002 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,771.098 ns |   678.6421 ns | 37.1987 ns | 64.95 |    0.86 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    42.664 ns |     5.7515 ns |  0.3153 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,020.153 ns |   218.3948 ns | 11.9710 ns | 47.35 |    0.39 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,957.291 ns | 1,073.6282 ns | 58.8492 ns | 69.32 |    1.27 | 0.1640 |    2776 B |          NA |
