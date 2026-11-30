```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.99GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  54.40 ns | 42.058 ns | 2.305 ns |  0.28 |      - |         - |        0.00 |
| ExistsAsync_True   |  62.77 ns |  1.525 ns | 0.084 ns |  0.32 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 196.45 ns | 17.840 ns | 0.978 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss | 131.10 ns |  3.680 ns | 0.202 ns |  0.67 |      - |         - |        0.00 |
