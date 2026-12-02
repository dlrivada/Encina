```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.47GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.1 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                         | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Policy: create (fast path)&#39;                   | 1,271.7 ns |   688.8 ns | 37.75 ns |  1.00 |    0.00 |    3 | 0.0744 | 0.0362 |    1248 B |        1.00 |
| &#39;Policy: get retention period (cached lookup)&#39; |   684.9 ns |   308.0 ns | 16.88 ns |  0.54 |    0.02 |    1 | 0.0391 | 0.0191 |     672 B |        0.54 |
| &#39;Policy: get by ID&#39;                            |   994.4 ns | 1,009.5 ns | 55.33 ns |  0.78 |    0.04 |    2 | 0.0515 | 0.0248 |     864 B |        0.69 |
| &#39;Policy: deactivate&#39;                           |   877.2 ns |   491.8 ns | 26.96 ns |  0.69 |    0.03 |    2 | 0.0401 | 0.0200 |     696 B |        0.56 |
