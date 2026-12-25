```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                         | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1.752 μs | 0.1137 μs | 0.1702 μs |  1.00 |    0.00 |    4 | 0.0725 | 0.0362 |    1248 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; | 1.009 μs | 0.0247 μs | 0.0361 μs |  0.58 |    0.06 |    1 | 0.0372 | 0.0191 |     640 B |        0.51 |
| &#39;Policy: get by ID&#39;                            | 1.351 μs | 0.0445 μs | 0.0666 μs |  0.78 |    0.08 |    3 | 0.0496 | 0.0248 |     864 B |        0.69 |
| &#39;Policy: deactivate&#39;                           | 1.164 μs | 0.0302 μs | 0.0452 μs |  0.67 |    0.06 |    2 | 0.0381 | 0.0191 |     680 B |        0.54 |
