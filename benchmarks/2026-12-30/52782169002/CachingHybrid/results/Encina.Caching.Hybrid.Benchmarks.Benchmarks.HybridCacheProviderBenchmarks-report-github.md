```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   893.3 ns |  53.12 ns | 2.91 ns |  0.83 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   968.3 ns |  92.43 ns | 5.07 ns |  0.90 | 0.0057 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,071.5 ns | 137.31 ns | 7.53 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   906.8 ns |  23.33 ns | 1.28 ns |  0.85 | 0.0067 |     624 B |        1.24 |
