```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  45.94 ns |  2.473 ns | 0.136 ns |  0.34 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.04 ns |  3.056 ns | 0.168 ns |  0.38 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 134.41 ns |  9.878 ns | 0.541 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 101.74 ns | 24.230 ns | 1.328 ns |  0.76 |      - |         - |        0.00 |
