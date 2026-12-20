```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |  35.25 ns | 0.329 ns | 0.493 ns |  0.33 |    0.01 |      - |         - |        0.00 |
| ExistsAsync_True   |  40.46 ns | 0.549 ns | 0.821 ns |  0.38 |    0.01 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 106.88 ns | 1.225 ns | 1.756 ns |  1.00 |    0.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  73.74 ns | 1.008 ns | 1.477 ns |  0.69 |    0.02 |      - |         - |        0.00 |
