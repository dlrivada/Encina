```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error          | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|---------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    26.4015 ns |      4.5153 ns |     0.2475 ns |  0.82 |    0.01 |      - |         - |          NA |
| TypeCheck_Cached               |     9.3995 ns |      1.9872 ns |     0.1089 ns |  0.29 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9564 ns |      0.0391 ns |     0.0021 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,031.8304 ns |    103.1879 ns |     5.6561 ns | 62.74 |    0.42 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    32.3844 ns |      4.2721 ns |     0.2342 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,419.9364 ns |    599.9229 ns |    32.8838 ns | 43.85 |    0.92 | 0.1316 |    2224 B |          NA |
| Send_Query_CacheHit            | 3,091.4112 ns | 21,203.1649 ns | 1,162.2170 ns | 95.46 |   31.09 | 0.1640 |    2776 B |          NA |
