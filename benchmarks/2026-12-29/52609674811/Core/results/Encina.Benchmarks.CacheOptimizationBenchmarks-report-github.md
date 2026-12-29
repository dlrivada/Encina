```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    34.125 ns |   2.1048 ns |  0.1154 ns |  0.80 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    11.607 ns |   2.5246 ns |  0.1384 ns |  0.27 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.127 ns |   0.0355 ns |  0.0019 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,532.558 ns | 414.8768 ns | 22.7408 ns | 59.16 |    0.55 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    42.807 ns |   4.6980 ns |  0.2575 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,991.190 ns | 306.0450 ns | 16.7754 ns | 46.52 |    0.42 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,708.218 ns | 710.4158 ns | 38.9403 ns | 63.27 |    0.85 | 0.1564 |    2680 B |          NA |
