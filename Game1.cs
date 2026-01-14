using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace johnnys_ship;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private int selectedCircleIndex = -1;

    private struct Circle
    {
        public Vector2 Center;
        public float Radius;
    }

    private Circle[] circles = new Circle[5];

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;

        _graphics.PreferredBackBufferWidth = 1000;
        _graphics.PreferredBackBufferHeight = 600;
    }

    private Circle ComputePentagonCenter(Vector2 A, Vector2 B, Vector2 C)
    {
        // Midpoints
        Vector2 midAC = (A + C) * 0.5f;
        Vector2 midAB = (A + B) * 0.5f;

        // Direction vectors
        Vector2 dirAC = C - A;
        Vector2 dirAB = B - A;

        // Perpendicular directions
        Vector2 perpAC = new Vector2(-dirAC.Y, dirAC.X);
        Vector2 perpAB = new Vector2(-dirAB.Y, dirAB.X);

        // Solve intersection of:
        // midAC + t * perpAC = midAB + u * perpAB
        float denominator = perpAC.X * perpAB.Y - perpAC.Y * perpAB.X;

        if (Math.Abs(denominator) < 1e-6f)
            throw new InvalidOperationException("Points are collinear or invalid for a regular pentagon.");

        Vector2 delta = midAB - midAC;

        float t = (delta.X * perpAB.Y - delta.Y * perpAB.X) / denominator;

        Vector2 center = midAC + t * perpAC;
        float radius = Vector2.Distance(center, A);

        return new Circle
        {
            Center = center,
            Radius = radius
        };
    }

    private void MakePentagon()
    {
        var pentagon = new Vector2[5] {
            new Vector2(0.0f,  1.0f),
            new Vector2(0.9510565f,  0.3090169f),
            new Vector2(0.5877852f, -0.8090169f),
            new Vector2(-0.5877852f, -0.8090169f),
            new Vector2(-0.9510565f,  0.3090169f)
        };

        for (int i = 0; i < 5; i++)
        {
            var point = pentagon[i] * 150 + Vector2.One * 400 - Vector2.UnitY * 50;

            circles[i] = new()
            {
                Center = point,
                Radius = 20
            };
        }
    }

    private void RandomizeCircles()
    {
        for (int i = 0; i < 5; i++)
        {
            circles[i] = new()
            {
                Center = new Vector2((float)Random.Shared.NextDouble() * 700 + 100, (float)Random.Shared.NextDouble() * 300 + 100),
                Radius = (float)Random.Shared.NextDouble() * 90 + 10
            };
        }
    }

    protected override void Initialize()
    {
        RandomizeCircles();

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        // TODO: use this.Content to load your game content here
    }

    protected override void Update(GameTime gameTime)
    {
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        if (Keyboard.GetState().IsKeyDown(Keys.A))
        {
            RandomizeCircles();
        }

        if (Keyboard.GetState().IsKeyDown(Keys.S))
        {
            MakePentagon();
        }

        var mouseState = Mouse.GetState();

        if (Keyboard.GetState().IsKeyDown(Keys.D))
        {
            var closestIndex = -1;
            var closestDistance = float.PositiveInfinity;
            var mousePoint = mouseState.Position;
            var mousePos = new Vector2(mousePoint.X, mousePoint.Y);

            for (int i = 0; i < 5; i++)
            {
                var circle = circles[i];
                var dist = Vector2.Distance(mousePos, circle.Center);

                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closestIndex = i;
                }
            }

            selectedCircleIndex = closestIndex;
        }

        if (mouseState.LeftButton == ButtonState.Pressed)
        {
            int targetIndex = 0;

            if (selectedCircleIndex >= 0)
            {
                targetIndex = selectedCircleIndex;
            }

            var circle = circles[targetIndex];
            var mousePos = mouseState.Position;
            circle.Center = new Vector2(mousePos.X, mousePos.Y);
            circles[targetIndex] = circle;
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);
        _spriteBatch.Begin();

        var furthestCenterDistance = 0f;
        var furthestDistance = 0f;
        Circle? furthestCircleA = null;
        var furthestCirclesFromA = new List<Circle>();

        for (int i = 0; i < 5; i++)
        {
            var circle = circles[i];
            LineUtility.DrawCircle(_spriteBatch, circle.Center, circle.Radius, Color.White, 2, 24);

            foreach (var refCircle in circles)
            {
                if (circle.Equals(refCircle)) continue;

                var centerDist = Vector2.Distance(circle.Center, refCircle.Center);
                var dist = centerDist - circle.Radius - refCircle.Radius;

                if (dist - furthestDistance > -0.01f)
                {
                    if (!circle.Equals(furthestCircleA))
                    {
                        furthestCircleA = circle;
                        furthestCirclesFromA.Clear();
                    }

                    furthestCirclesFromA.Add(refCircle);
                    furthestCenterDistance = centerDist;
                    furthestDistance = dist;
                }
            }
        }

        var circleA = (Circle)furthestCircleA;
        Vector2 shipPos;

        if (furthestCirclesFromA.Count == 1)
        {
            var furthestCircle = furthestCirclesFromA[0];
            var diffToFurthest = furthestCircle.Center - circleA.Center;
            var dirToFurthest = diffToFurthest;
            dirToFurthest.Normalize();
            var circleAEdge = circleA.Center + dirToFurthest * circleA.Radius;
            var furthestEdge = furthestCircle.Center - dirToFurthest * furthestCircle.Radius;

            shipPos = (circleAEdge + furthestEdge) / 2;
        }
        else
        {
            var furthestOne = furthestCirclesFromA[0];
            var furthestTwo = furthestCirclesFromA[1];
            shipPos = ComputePentagonCenter(circleA.Center, furthestOne.Center, furthestTwo.Center).Center;
        }

        var markerSize = 10;
        LineUtility.DrawLine(_spriteBatch, shipPos + new Vector2(0, -markerSize), shipPos + new Vector2(0, markerSize), Color.Red, 2);
        LineUtility.DrawLine(_spriteBatch, shipPos + new Vector2(-markerSize, 0), shipPos + new Vector2(markerSize, 0), Color.Red, 2);

        // total circle center average for reference
        var totalSumPos = Vector2.Zero;

        foreach (var circle in circles)
        {
            totalSumPos += circle.Center;
        }

        var avgTotalCenter = totalSumPos / 5;

        LineUtility.DrawLine(_spriteBatch, avgTotalCenter + new Vector2(-markerSize), avgTotalCenter + new Vector2(markerSize), Color.Orange, 2);
        LineUtility.DrawLine(_spriteBatch, avgTotalCenter + new Vector2(-markerSize, markerSize), avgTotalCenter + new Vector2(markerSize, -markerSize), Color.Orange, 2);

        // Dot32's solution
        Vector2 point = avgTotalCenter;
        for (int i = 0; i < 96; i++)
        {
            double value = FunctionAtPoint(point);
            double valuePlusX = FunctionAtPoint(new Vector2(point.X + 1.0f, point.Y));
            double valuePlusY = FunctionAtPoint(new Vector2(point.X, point.Y + 1.0f));
            float xDiff = (float)(value - valuePlusX);
            float yDiff = (float)(value - valuePlusY);
            float movement = 10;
            if (i > 16) {
                movement = 5;
            } else if (i > 32) {
                movement = 3;
            } else if (i > 50) {
                movement = 1;
            }
            point += new Vector2(xDiff * movement, yDiff * movement);

            // Debug intermediate steps
            if (i % 8 == 0) {
                LineUtility.DrawLine(_spriteBatch, point + new Vector2(0, -markerSize), point + new Vector2(0, markerSize), Color.Green, 2);
                LineUtility.DrawLine(_spriteBatch, point + new Vector2(-markerSize, 0), point + new Vector2(markerSize, 0), Color.Green, 2);
            }
        }

        LineUtility.DrawLine(_spriteBatch, point + new Vector2(-markerSize), point + new Vector2(markerSize), Color.White, 2);
        LineUtility.DrawLine(_spriteBatch, point + new Vector2(-markerSize, markerSize), point + new Vector2(markerSize, -markerSize), Color.White, 2);

        _spriteBatch.End();

        base.Draw(gameTime);
    }

    private double FunctionAtPoint(Vector2 p) {
        double distance = 0;
        foreach (var circle in circles) 
        {
            double current = SdCircle(- circle.Center + p, circle.Radius);
            distance = Math.Max(distance, current);
        }
        return distance;
    }

    private double SdCircle(Vector2 p, double r) {
        return p.Length() - r;
    }
}