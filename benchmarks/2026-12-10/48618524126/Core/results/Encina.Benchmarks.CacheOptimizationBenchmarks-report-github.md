```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    26.4287 ns |  11.3400 ns |  0.6216 ns |  0.84 |    0.02 |      - |         - |          NA |
| TypeCheck_Cached               |     9.6296 ns |   0.7000 ns |  0.0384 ns |  0.31 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9687 ns |   0.0886 ns |  0.0049 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,990.3496 ns | 133.8920 ns |  7.3391 ns | 63.40 |    1.24 | 0.1602 |    2704 B |          NA |
| Cache_GetOrAdd_Direct          |    31.4030 ns |  12.8327 ns |  0.7034 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,460.0231 ns | 487.2876 ns | 26.7099 ns | 46.51 |    1.16 | 0.1221 |    2064 B |          NA |
| Send_Query_CacheHit            | 2,113.9416 ns | 319.7766 ns | 17.5280 ns | 67.34 |    1.39 | 0.1564 |    2680 B |          NA |
