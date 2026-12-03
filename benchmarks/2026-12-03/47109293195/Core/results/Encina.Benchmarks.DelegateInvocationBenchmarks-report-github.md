```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error       | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|------------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     30.36 ns |    11.03 ns |   0.605 ns |     1.34 |    0.06 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     22.71 ns |    22.24 ns |   1.219 ns |     1.00 |    0.00 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 55,943.90 ns | 3,512.12 ns | 192.511 ns | 2,468.22 |  111.81 | 0.3052 | 0.2441 |    5287 B |       47.21 |
| GenericTypeConstruction |    103.49 ns |    40.17 ns |   2.202 ns |     4.57 |    0.22 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     67.10 ns |    13.72 ns |   0.752 ns |     2.96 |    0.14 | 0.0105 |      - |     176 B |        1.57 |
