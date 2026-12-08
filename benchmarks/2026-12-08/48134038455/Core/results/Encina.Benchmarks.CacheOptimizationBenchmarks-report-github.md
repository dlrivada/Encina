```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    35.482 ns |   2.0687 ns |  0.1134 ns |  0.82 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    12.026 ns |   1.2784 ns |  0.0701 ns |  0.28 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.144 ns |   0.0172 ns |  0.0009 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,762.149 ns |  75.0765 ns |  4.1152 ns | 63.65 |    0.30 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    43.396 ns |   4.1013 ns |  0.2248 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,027.161 ns | 248.5029 ns | 13.6213 ns | 46.71 |    0.34 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,900.853 ns | 315.9272 ns | 17.3170 ns | 66.85 |    0.46 | 0.1640 |    2776 B |          NA |
