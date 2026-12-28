```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.71 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   997.6 ns | 155.72 ns |  8.54 ns |  0.82 | 0.0057 |     624 B |        1.24 |
| ExistsAsync_True   | 1,051.5 ns |  70.62 ns |  3.87 ns |  0.86 | 0.0057 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,222.7 ns |  59.87 ns |  3.28 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1,026.4 ns | 228.98 ns | 12.55 ns |  0.84 | 0.0057 |     624 B |        1.24 |
