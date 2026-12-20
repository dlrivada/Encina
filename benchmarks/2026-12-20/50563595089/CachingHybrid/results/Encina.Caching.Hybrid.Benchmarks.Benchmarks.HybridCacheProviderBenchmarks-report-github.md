```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean       | Error   | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|--------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   904.9 ns | 4.39 ns |  6.44 ns |  0.85 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   944.6 ns | 9.70 ns | 14.52 ns |  0.89 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,067.3 ns | 4.88 ns |  6.68 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   932.9 ns | 4.29 ns |  6.42 ns |  0.87 | 0.0067 |     624 B |        1.24 |
