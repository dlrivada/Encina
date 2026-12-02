```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean          | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |--------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    27.3807 ns |    10.6091 ns |  0.5815 ns |  0.87 |    0.02 |      - |         - |          NA |
| TypeCheck_Cached               |     9.4713 ns |     1.6241 ns |  0.0890 ns |  0.30 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     0.9372 ns |     0.6820 ns |  0.0374 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 1,977.3399 ns |   147.8327 ns |  8.1032 ns | 63.01 |    1.06 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    31.3897 ns |    10.9927 ns |  0.6025 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 1,405.4573 ns |   345.9816 ns | 18.9644 ns | 44.79 |    0.90 | 0.1316 |    2224 B |          NA |
| Send_Query_CacheHit            | 2,163.5134 ns | 1,219.5263 ns | 66.8464 ns | 68.94 |    2.17 | 0.1640 |    2776 B |          NA |
