```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean      | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |  53.65 ns |  2.384 ns | 0.131 ns |  0.29 |      - |         - |        0.00 |
| ExistsAsync_True   |  66.51 ns |  1.250 ns | 0.068 ns |  0.35 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 187.95 ns | 20.113 ns | 1.102 ns |  1.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 129.72 ns |  4.763 ns | 0.261 ns |  0.69 |      - |         - |        0.00 |
