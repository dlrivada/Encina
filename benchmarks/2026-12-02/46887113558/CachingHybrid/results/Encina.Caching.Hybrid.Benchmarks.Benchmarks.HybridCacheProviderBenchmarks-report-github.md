```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.7 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   909.4 ns |  71.47 ns | 3.92 ns |  0.83 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   941.2 ns |  39.39 ns | 2.16 ns |  0.86 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,095.9 ns | 107.24 ns | 5.88 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   902.5 ns |  74.59 ns | 4.09 ns |  0.82 | 0.0067 |     624 B |        1.24 |
