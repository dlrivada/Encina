```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.38 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                               | Mean       | Error    | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------- |-----------:|---------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Record: track entity&#39;               | 1,604.9 ns | 46.98 ns | 70.32 ns |  1.00 |    0.00 |    2 | 0.0114 | 0.0095 |    1088 B |        1.00 |
| &#39;Record: mark expired&#39;               |   996.1 ns | 19.41 ns | 27.84 ns |  0.62 |    0.03 |    1 | 0.0057 | 0.0038 |     608 B |        0.56 |
| &#39;Record: mark deleted (terminal)&#39;    | 1,012.5 ns | 56.51 ns | 82.83 ns |  0.63 |    0.06 |    1 | 0.0067 | 0.0057 |     592 B |        0.54 |
| &#39;Record: mark anonymized (terminal)&#39; | 1,045.7 ns | 24.92 ns | 37.30 ns |  0.65 |    0.04 |    1 | 0.0067 | 0.0057 |     592 B |        0.54 |
