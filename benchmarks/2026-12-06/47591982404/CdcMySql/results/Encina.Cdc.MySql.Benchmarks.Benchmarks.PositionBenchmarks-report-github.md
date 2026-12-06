```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|-----------:|------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.953 ns |  0.0212 ns |  0.0298 ns |  0.59 |    0.05 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.699 ns |  0.3752 ns |  0.5499 ns |  1.00 |    0.00 | 0.0005 |      40 B |        1.00 |
| FromBytes            | 548.342 ns | 14.0078 ns | 19.6369 ns | 82.36 |    6.98 | 0.0076 |     688 B |       17.20 |
| ToBytes              | 636.090 ns |  7.6867 ns | 10.5217 ns | 95.54 |    7.53 | 0.0057 |     504 B |       12.60 |
