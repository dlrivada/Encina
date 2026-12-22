```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.21 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.81 ns | 10.652 ns | 0.584 ns |  0.31 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.97 ns |  4.790 ns | 0.263 ns |  0.36 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 142.62 ns | 55.170 ns | 3.024 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 101.33 ns | 21.331 ns | 1.169 ns |  0.71 |      - |         - |        0.00 |
