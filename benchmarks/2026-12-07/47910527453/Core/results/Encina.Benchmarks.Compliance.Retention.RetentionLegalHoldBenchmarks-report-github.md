```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.19GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error      | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|-----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1,239.9 ns |   653.6 ns | 35.83 ns |  1.00 |    0.00 |    2 | 0.0114 | 0.0095 |     960 B |        1.00 |
| &#39;Legal hold: lift&#39;                         |   978.2 ns | 1,142.2 ns | 62.61 ns |  0.79 |    0.05 |    1 | 0.0076 | 0.0067 |     696 B |        0.72 |
| &#39;Legal hold: has active holds (read-only)&#39; |   841.7 ns |   913.1 ns | 50.05 ns |  0.68 |    0.04 |    1 | 0.0067 | 0.0057 |     592 B |        0.62 |
