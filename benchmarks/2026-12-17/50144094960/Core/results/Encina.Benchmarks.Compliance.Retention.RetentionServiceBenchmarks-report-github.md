```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.34 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,648.3 ns |   733.1 ns | 40.19 ns |  1.00 |    0.00 |    3 | 0.0134 | 0.0114 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   902.4 ns |   409.6 ns | 22.45 ns |  0.55 |    0.02 |    1 | 0.0067 | 0.0057 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            | 1,379.8 ns | 1,494.9 ns | 81.94 ns |  0.84 |    0.05 |    2 | 0.0095 | 0.0076 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1,048.4 ns |   669.4 ns | 36.69 ns |  0.64 |    0.02 |    1 | 0.0076 | 0.0057 |     648 B |        0.53 |
