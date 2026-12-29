```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                                     | Mean       | Error     | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |-----------:|----------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1,538.6 ns | 625.11 ns | 34.26 ns |  1.00 |    0.00 |    3 | 0.0095 | 0.0076 |     928 B |        1.00 |
| &#39;Legal hold: lift&#39;                         | 1,180.1 ns | 207.66 ns | 11.38 ns |  0.77 |    0.02 |    2 | 0.0076 | 0.0057 |     648 B |        0.70 |
| &#39;Legal hold: has active holds (read-only)&#39; |   962.1 ns |  17.60 ns |  0.96 ns |  0.63 |    0.01 |    1 | 0.0057 | 0.0048 |     560 B |        0.60 |
