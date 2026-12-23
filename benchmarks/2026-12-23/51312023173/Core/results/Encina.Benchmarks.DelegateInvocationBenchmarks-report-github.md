```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.62 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|----------:|------------:|
| CompiledDelegate        |     31.30 ns |     6.742 ns |   0.370 ns |     1.87 |    0.02 | 0.0010 |      80 B |        1.00 |
| DirectCall              |     16.77 ns |     0.543 ns |   0.030 ns |     1.00 |    0.00 | 0.0009 |      80 B |        1.00 |
| ExpressionCompilation   | 34,525.29 ns | 3,720.852 ns | 203.952 ns | 2,058.24 |   11.00 | 0.0610 |    5287 B |       66.09 |
| GenericTypeConstruction |    116.93 ns |    12.259 ns |   0.672 ns |     6.97 |    0.04 | 0.0017 |     144 B |        1.80 |
| MethodInfoInvoke        |     75.57 ns |     1.917 ns |   0.105 ns |     4.51 |    0.01 | 0.0017 |     144 B |        1.80 |
