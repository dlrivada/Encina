```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.6 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.356 ns |  0.1421 ns | 0.0078 ns |  0.52 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   8.352 ns |  1.1154 ns | 0.0611 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 581.094 ns |  7.8336 ns | 0.4294 ns | 69.58 |    0.44 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 682.325 ns | 50.7781 ns | 2.7833 ns | 81.70 |    0.59 | 0.0057 |     504 B |       12.60 |
