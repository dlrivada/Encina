```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev    | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|----------:|---------:|--------:|-------:|----------:|------------:|
| CompiledDelegate        |     31.62 ns |     3.847 ns |  0.211 ns |     1.65 |    0.01 | 0.0010 |      80 B |        1.00 |
| DirectCall              |     19.16 ns |     0.890 ns |  0.049 ns |     1.00 |    0.00 | 0.0009 |      80 B |        1.00 |
| ExpressionCompilation   | 34,388.49 ns | 1,682.839 ns | 92.242 ns | 1,794.50 |    5.75 | 0.0610 |    5287 B |       66.09 |
| GenericTypeConstruction |    122.13 ns |    13.109 ns |  0.719 ns |     6.37 |    0.04 | 0.0017 |     144 B |        1.80 |
| MethodInfoInvoke        |     81.07 ns |     6.638 ns |  0.364 ns |     4.23 |    0.02 | 0.0017 |     144 B |        1.80 |
