```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.07GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.15 ns |  0.464 ns | 0.025 ns |  0.31 |      - |         - |        0.00 |
| ExistsAsync_True   |  48.93 ns |  0.974 ns | 0.053 ns |  0.35 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 140.96 ns | 16.309 ns | 0.894 ns |  1.00 | 0.0017 |     144 B |        1.00 |
| GetAsync_CacheMiss |  93.08 ns |  1.935 ns | 0.106 ns |  0.66 |      - |         - |        0.00 |
