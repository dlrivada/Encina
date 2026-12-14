```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.75 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error      | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|-----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |   851.3 ns |   440.3 ns | 24.13 ns |  0.85 |    0.02 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   893.5 ns |   665.8 ns | 36.49 ns |  0.89 |    0.03 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,002.1 ns |   207.8 ns | 11.39 ns |  1.00 |    0.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   891.1 ns | 1,027.2 ns | 56.30 ns |  0.89 |    0.05 | 0.0067 |     624 B |        1.24 |
