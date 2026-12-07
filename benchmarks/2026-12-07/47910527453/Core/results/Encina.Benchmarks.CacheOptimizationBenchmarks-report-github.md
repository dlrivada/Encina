```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.11 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error       | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    33.6623 ns |   0.7616 ns |  0.0417 ns |  0.83 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    11.9633 ns |   0.0722 ns |  0.0040 ns |  0.29 |    0.00 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9327 ns |   0.0586 ns |  0.0032 ns |  0.02 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,303.4958 ns | 218.8710 ns | 11.9971 ns | 56.68 |    0.27 | 0.0305 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    40.6387 ns |   1.3174 ns |  0.0722 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,606.5481 ns | 114.0826 ns |  6.2533 ns | 39.53 |    0.15 | 0.0248 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,392.6747 ns |  36.7376 ns |  2.0137 ns | 58.88 |    0.10 | 0.0305 |    2776 B |          NA |
