```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.29 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                         | Mean         | Error         | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |-------------:|--------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Cache_TryGetValue_ThenGetOrAdd |    34.166 ns |     1.6990 ns |  0.0931 ns |  0.78 |    0.00 |      - |         - |          NA |
| TypeCheck_Cached               |    12.228 ns |     5.1415 ns |  0.2818 ns |  0.28 |    0.01 |      - |         - |          NA |
| TypeCheck_Direct               |     1.144 ns |     0.0299 ns |  0.0016 ns |  0.03 |    0.00 |      - |         - |          NA |
| Send_Command_CacheHit          | 2,974.230 ns | 1,232.0490 ns | 67.5328 ns | 68.33 |    1.37 | 0.1640 |    2800 B |          NA |
| Cache_GetOrAdd_Direct          |    43.528 ns |     3.7081 ns |  0.2033 ns |  1.00 |    0.00 |      - |         - |          NA |
| Publish_Notification_CacheHit  | 2,118.593 ns |   192.4099 ns | 10.5466 ns | 48.67 |    0.29 | 0.1297 |    2224 B |          NA |
| Send_Query_CacheHit            | 3,073.023 ns |   193.9776 ns | 10.6326 ns | 70.60 |    0.36 | 0.1640 |    2776 B |          NA |
