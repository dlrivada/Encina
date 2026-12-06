```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.37 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                     | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Legal hold: place (cross-aggregate)&#39;      | 1.644 μs | 0.0208 μs | 0.0312 μs |  1.00 |    0.00 |    3 | 0.0114 | 0.0095 |     992 B |        1.00 |
| &#39;Legal hold: lift&#39;                         | 1.186 μs | 0.0148 μs | 0.0222 μs |  0.72 |    0.02 |    2 | 0.0076 | 0.0057 |     712 B |        0.72 |
| &#39;Legal hold: has active holds (read-only)&#39; | 1.006 μs | 0.0085 μs | 0.0121 μs |  0.61 |    0.01 |    1 | 0.0067 | 0.0057 |     592 B |        0.60 |
