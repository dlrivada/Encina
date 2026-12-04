```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.78GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.36 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    46.548 ns |     5.0038 ns |  0.2743 ns |  0.84 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.265 ns |     1.8681 ns |  0.1024 ns |  0.28 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.452 ns |     0.0288 ns |  0.0016 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,653.809 ns | 1,133.7910 ns | 62.1469 ns | 65.86 |    1.07 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    55.482 ns |     8.1125 ns |  0.4447 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,635.592 ns |   471.4710 ns | 25.8429 ns | 47.51 |    0.52 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 3,756.138 ns |   127.7003 ns |  6.9997 ns | 67.70 |    0.48 | 0.1602 |    2776 B |          NA |
