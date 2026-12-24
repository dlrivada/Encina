```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error    | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|---------:|--------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   912.3 ns |  7.46 ns | 0.41 ns |  0.84 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   931.1 ns | 62.86 ns | 3.45 ns |  0.86 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,081.6 ns | 54.27 ns | 2.97 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   903.1 ns | 21.10 ns | 1.16 ns |  0.83 | 0.0067 |     624 B |        1.24 |
