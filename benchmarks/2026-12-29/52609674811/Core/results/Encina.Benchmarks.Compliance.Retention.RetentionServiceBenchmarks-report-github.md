```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.51 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,848.7 ns | 2,360.0 ns | 129.36 ns |  1.00 |    0.00 |    4 | 0.0725 | 0.0343 |    1216 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   948.8 ns |   464.6 ns |  25.46 ns |  0.51 |    0.03 |    1 | 0.0372 | 0.0191 |     640 B |        0.53 |
| &#39;Policy: get by ID&#39;                            | 1,399.6 ns |   786.6 ns |  43.11 ns |  0.76 |    0.05 |    3 | 0.0496 | 0.0248 |     832 B |        0.68 |
| &#39;Policy: deactivate&#39;                           | 1,144.6 ns |   191.4 ns |  10.49 ns |  0.62 |    0.04 |    2 | 0.0381 | 0.0191 |     648 B |        0.53 |
