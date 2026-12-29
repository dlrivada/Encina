```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.49 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error        | StdDev     | Ratio    | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-------------:|-----------:|---------:|--------:|-------:|----------:|------------:|
| CompiledDelegate        |     30.31 ns |     7.674 ns |   0.421 ns |     1.60 |    0.02 | 0.0032 |      80 B |        1.00 |
| DirectCall              |     18.95 ns |     2.613 ns |   0.143 ns |     1.00 |    0.00 | 0.0032 |      80 B |        1.00 |
| ExpressionCompilation   | 65,880.63 ns | 2,439.532 ns | 133.719 ns | 3,477.40 |   23.54 | 0.1221 |    5270 B |       65.88 |
| GenericTypeConstruction |    115.24 ns |     0.884 ns |   0.048 ns |     6.08 |    0.04 | 0.0057 |     144 B |        1.80 |
| MethodInfoInvoke        |     75.38 ns |     1.887 ns |   0.103 ns |     3.98 |    0.03 | 0.0057 |     144 B |        1.80 |
