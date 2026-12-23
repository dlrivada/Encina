```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   894.3 ns |  52.02 ns |  2.85 ns |  0.82 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   945.8 ns |  47.57 ns |  2.61 ns |  0.86 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,094.4 ns | 266.53 ns | 14.61 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   905.9 ns |  35.98 ns |  1.97 ns |  0.83 | 0.0067 |     624 B |        1.24 |
