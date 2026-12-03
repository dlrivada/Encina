```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|------------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,589.1 ns | 1,502.47 ns | 82.36 ns |  1.00 |    0.00 |    3 | 0.0134 | 0.0114 |    1248 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   884.6 ns |   423.60 ns | 23.22 ns |  0.56 |    0.03 |    1 | 0.0076 | 0.0067 |     672 B |        0.54 |
| &#39;Policy: get by ID&#39;                            | 1,173.5 ns |    88.42 ns |  4.85 ns |  0.74 |    0.03 |    2 | 0.0095 | 0.0076 |     864 B |        0.69 |
| &#39;Policy: deactivate&#39;                           |   955.0 ns | 1,386.86 ns | 76.02 ns |  0.60 |    0.05 |    1 | 0.0076 | 0.0057 |     680 B |        0.54 |
