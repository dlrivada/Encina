```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                         | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,579.6 ns | 56.99 ns | 85.30 ns |  1.00 |    0.00 |    4 | 0.0744 | 0.0362 |    1280 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   742.9 ns | 37.22 ns | 54.56 ns |  0.47 |    0.04 |    1 | 0.0391 | 0.0191 |     672 B |        0.53 |
| &#39;Policy: get by ID&#39;                            | 1,150.0 ns | 51.12 ns | 76.51 ns |  0.73 |    0.06 |    3 | 0.0515 | 0.0248 |     896 B |        0.70 |
| &#39;Policy: deactivate&#39;                           |   971.5 ns | 45.12 ns | 66.14 ns |  0.62 |    0.05 |    2 | 0.0401 | 0.0200 |     696 B |        0.54 |
