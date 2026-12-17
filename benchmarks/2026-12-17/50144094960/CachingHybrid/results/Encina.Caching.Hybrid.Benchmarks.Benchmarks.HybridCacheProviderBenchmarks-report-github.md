```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |   878.7 ns | 818.24 ns | 44.85 ns |  0.78 |    0.04 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   883.3 ns |  19.49 ns |  1.07 ns |  0.78 |    0.02 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,133.8 ns | 645.80 ns | 35.40 ns |  1.00 |    0.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   851.0 ns |   1.78 ns |  0.10 ns |  0.75 |    0.02 | 0.0067 |     624 B |        1.24 |
