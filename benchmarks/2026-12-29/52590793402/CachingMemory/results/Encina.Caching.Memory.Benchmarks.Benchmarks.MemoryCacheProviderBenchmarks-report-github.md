```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  47.04 ns |  2.820 ns | 0.155 ns |  0.32 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.33 ns |  2.628 ns | 0.144 ns |  0.35 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 144.83 ns | 12.401 ns | 0.680 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  99.15 ns |  1.340 ns | 0.073 ns |  0.68 |      - |         - |        0.00 |
