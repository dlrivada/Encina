```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.05GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.31 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    43.488 ns |   1.0047 ns |  0.0551 ns |  0.84 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    15.068 ns |   1.2774 ns |  0.0700 ns |  0.29 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.305 ns |   0.0719 ns |  0.0039 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,837.565 ns | 591.4791 ns | 32.4210 ns | 74.13 |    0.69 | 0.1602 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    51.772 ns |   6.1782 ns |  0.3386 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,663.381 ns | 140.4040 ns |  7.6960 ns | 51.45 |    0.32 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 3,925.987 ns |  52.4110 ns |  2.8728 ns | 75.83 |    0.43 | 0.1602 |    2776 B |          NA |
