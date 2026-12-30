```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.557 ns |  0.2544 ns | 0.0139 ns |  0.56 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |   8.120 ns |  4.8375 ns | 0.2652 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 580.402 ns | 20.7673 ns | 1.1383 ns | 71.53 |    2.03 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 672.807 ns | 27.9528 ns | 1.5322 ns | 82.92 |    2.35 | 0.0057 |     504 B |       12.60 |
