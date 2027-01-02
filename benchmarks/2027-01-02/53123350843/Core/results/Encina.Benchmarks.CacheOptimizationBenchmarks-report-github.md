```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    41.486 ns |   9.0411 ns |  0.4956 ns |  0.85 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |    15.472 ns |   2.5266 ns |  0.1385 ns |  0.32 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     1.304 ns |   0.0012 ns |  0.0001 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 3,598.014 ns | 153.2716 ns |  8.4013 ns | 73.80 |    0.16 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    48.754 ns |   0.7468 ns |  0.0409 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,738.233 ns | 318.6563 ns | 17.4666 ns | 56.16 |    0.31 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 3,788.176 ns |  50.5025 ns |  2.7682 ns | 77.70 |    0.07 | 0.1564 |    2680 B |          NA |
