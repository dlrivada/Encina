```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.13 ns |  1.875 ns | 0.103 ns |  0.32 |      - |         - |        0.00 |
| ExistsAsync_True   |  48.81 ns |  1.549 ns | 0.085 ns |  0.35 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 137.94 ns | 17.590 ns | 0.964 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss |  93.10 ns |  3.380 ns | 0.185 ns |  0.67 |      - |         - |        0.00 |
