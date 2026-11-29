```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean     | Error    | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|---------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 33.86 ns | 0.050 ns | 0.070 ns |  0.34 |      - |         - |        0.00 |
| ExistsAsync_True   | 38.16 ns | 0.053 ns | 0.078 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 99.43 ns | 0.680 ns | 1.018 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 73.12 ns | 0.192 ns | 0.282 ns |  0.74 |      - |         - |        0.00 |
