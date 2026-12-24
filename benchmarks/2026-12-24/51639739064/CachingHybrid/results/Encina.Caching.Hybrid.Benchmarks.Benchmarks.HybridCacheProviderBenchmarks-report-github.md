```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|----------:|--------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  |   911.5 ns |  60.80 ns | 3.33 ns |  0.84 | 0.0067 |     624 B |        1.24 |
| ExistsAsync_True   |   938.0 ns |  26.53 ns | 1.45 ns |  0.87 | 0.0067 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,079.3 ns | 117.02 ns | 6.41 ns |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss |   902.8 ns |  39.54 ns | 2.17 ns |  0.84 | 0.0067 |     624 B |        1.24 |
